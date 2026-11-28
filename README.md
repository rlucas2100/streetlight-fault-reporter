# Report a streetlight fault

A council-style digital service built with **ASP.NET Core Razor Pages, EF Core and SQLite**.
Residents report a streetlight that is out, flickering or on during the day, and can mark it
on a map of Wandsworth and Richmond. The street lighting team triages the reports in a staff
queue and on a staff map, and other systems can use a small JSON and GeoJSON API.

> **This is a portfolio demo.** The reports, staff and phone number are fictional, and nothing
> is sent to a council. Street names and map positions are real places around Balham,
> Wandsworth and Richmond.

![The start page: a pixel art terrace at night where one streetlight is out and a resident is reporting it](docs/screenshots/start-page.png)

## What it does

| Screen | What happens |
| --- | --- |
| **Report a fault** | The resident gives the street and the nearest landmark, picks what is wrong (light out, flickering or on during daylight) and can add the lamp post number and a description. They can also drop a pin on a map, or use their location. |
| **Confirmation** | Shows a reference such as `SL-7K4M2Q`, the location they reported and their pin. |
| **Staff queue** | Signed-in staff filter reports by status, search by reference, street or landmark, and open a report. |
| **Staff map** | Every report with a pin, as traffic light coloured pixel art markers, plus a list of reports without one. |
| **Report detail** | Staff move a report from Received to In progress to Resolved, with an optional note. Every change is recorded with who made it and when. A mini map shows the pin. |
| **JSON API** | `GET /api/reports`, `GET /api/reports/{reference}`, `POST /api/reports` and a GeoJSON map layer at `/api/reports.geojson`, described by an OpenAPI document. |

<p>
  <img src="docs/screenshots/report-form.png" width="49%" alt="The report form with a map: the resident's pin on Balham High Road, a suggested street name, and a notice that a fault near here is already reported">
  <img src="docs/screenshots/confirmation.png" width="49%" alt="The confirmation page, showing the reference number in a large amber box and a mini map of the pin">
</p>
<p>
  <img src="docs/screenshots/staff-queue.png" width="49%" alt="The staff queue: a table of reports with traffic light status tags">
  <img src="docs/screenshots/staff-report.png" width="49%" alt="A report's detail page with a mini map, its history and a traffic light progress indicator">
</p>

![The staff map: pixel art pins across Balham, Wandsworth, Putney and Richmond, coloured red, amber and green by status](docs/screenshots/staff-map.png)

## Design decisions

- **The lamp post number is optional.** Someone standing on a dark street often cannot read the
  small plate on the post, so the form asks for a landmark instead ("outside the library,
  opposite the bus stop"). The number helps, but nobody is blocked without it.
- **The map is optional too.** Words are always enough. The map only appears once JavaScript is
  running, a single tap places the pin (nothing needs dragging), keyboard users get a crosshair
  and a "put the pin in the middle" button, and residents at the light can use their location.
- **Fewer duplicate reports.** When a pin lands within 80 metres of a fault that is already
  reported, the form says so, so residents know they need not report it again.
- **A suggested street name, done carefully.** The server asks OpenStreetMap's Nominatim service
  which street the pin is on. Answers are cached, and the whole app is limited to one lookup a
  second to respect Nominatim's usage policy. Only places in the service area are looked up, and
  if the lookup fails the form simply carries on without a suggestion.
- **References are random and easy to read aloud.** `SL-7K4M2Q` is generated with a
  cryptographic random number generator, so references cannot be guessed or worked through in
  order. It leaves out 0/O, 1/I/L and U, so it reads clearly over the phone and is unlikely to
  spell a word.
- **Statuses are a traffic light.** Red for Received, amber for In progress, green for Resolved.
  As on a real traffic light, the position of the lit lamp carries the meaning as well as the
  colour. Map pins carry a symbol (!, ... or a tick) as well as a colour, and the status is always
  written out in words.
- **No personal data.** The form never asks for a name or email address. Descriptions are kept
  out of the public API and out of the logs, in case residents type personal details into them.
- **Pixel art drawn as text.** The illustrations and map pins are ASCII art in
  [`SpriteLibrary.cs`](src/StreetlightReports/PixelArt/SpriteLibrary.cs), turned into inline SVG
  by a custom tag helper (`<pixel-sprite name="lamp-out" />`). They are sharp at any size, need
  no image files, and the stylesheet can animate or recolour parts of them.

## Accessibility (WCAG 2.2 AA)

Built to meet WCAG 2.2 at level AA, following patterns from the GOV.UK Design System.

| What | How |
| --- | --- |
| Forms | Visible labels, hints and errors linked with `aria-describedby`; an error summary that links to each field and lists every problem at once; "Error:" added to the page title; answers (including the pin) kept after a failed submit (3.3.7 Redundant Entry). |
| Maps | Optional, with a text alternative everywhere. Tap to place a pin instead of dragging (2.5.7 Dragging Movements); arrow keys, a crosshair and Enter for keyboard users; status messages read out by screen readers; pins differ by symbol as well as colour. |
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
| A01 Broken access control | The whole `/Staff` folder needs the Staff role. The confirmation page reads the reference from an encrypted cookie, not the URL. The street lookup only ever calls one fixed host, for points inside the service area, so it cannot be used for server-side request forgery. |
| A02 Security misconfiguration | Content Security Policy with no inline scripts or styles (images only from this site and OpenStreetMap's tile server), `nosniff`, `frame-ancestors 'none'`, HSTS, and no stack traces outside development. |
| A03 Software supply chain failures | Few dependencies, pinned versions, `dotnet list package --vulnerable` checks, and the font and Leaflet are hosted here rather than on a CDN. Leaflet's download was checked against the checksum published on npm. |
| A04 Cryptographic failures | HTTPS only. Passwords are salted and hashed by ASP.NET Core Identity. Cookies are encrypted with Data Protection. |
| A05 Injection | EF Core always sends values as SQL parameters, Razor encodes all output, map pop-ups are built with `textContent` rather than HTML strings, and the CSP blocks inline script. |
| A06 Insecure design | Rate limits on reports, sign-in and street lookups, a separate input model to stop over-posting, and checks that stop two staff members overwriting each other's changes. |
| A07 Authentication failures | Account lockout after 5 attempts, long passwords (NCSC guidance), one generic error message, `__Host-` cookies that are `Secure`, `HttpOnly` and `SameSite`, sign-out by POST only, and protection against open redirects. |
| A08 Software or data integrity failures | Anti-forgery tokens on every form, a database `CHECK` constraint so a pin is always complete, and a status history that is only ever appended to. |
| A09 Security logging and alerting failures | Failed sign-ins, status changes and failed street lookups are logged; personal data is not. |
| A10 Mishandling of exceptional conditions | Friendly error pages, JSON problem details for the API, status changes that fail closed when the data has moved on, and a street lookup that degrades gracefully when Nominatim is slow or down. |

## Tech stack

- **.NET 10** (long-term support): ASP.NET Core Razor Pages and minimal APIs
- **EF Core 10** with **SQLite** (one line to change for SQL Server)
- **ASP.NET Core Identity** for staff accounts
- **Leaflet 1.9** with **OpenStreetMap** tiles for maps, and **Nominatim** for street names
- **xUnit** and `WebApplicationFactory`: 73 unit and integration tests
- Hand-written CSS and a small amount of vanilla JavaScript for progressive enhancement. Every page works without JavaScript.

## Running it locally

You need the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```bash
git clone https://github.com/rlucas2100/streetlight-fault-reporter.git
cd streetlight-fault-reporter

# Trust the local HTTPS certificate (once per machine)
dotnet dev-certs https --trust

# Choose a password for the demo staff account. It is stored outside the repository.
dotnet user-secrets set "DemoStaff:Password" "choose-a-long-passphrase" --project src/StreetlightReports

dotnet run --project src/StreetlightReports
```

Open <https://localhost:7115>. To see the staff area, sign in as `staff@example.org` with the
password you chose.

The SQLite database is created and filled with fictional reports on first run, at
`src/StreetlightReports/App_Data/streetlights.db`. Delete that file to start again. If you ran
an earlier version, delete it once so the demo reports come back with their map pins.

## Running the tests

```bash
dotnet test
```

The integration tests start the real app in memory with a throwaway database. They cover the resident journey,
map pins, anti-forgery protection, over-posting, staff sign-in, the status rules, the API, the GeoJSON layer and
the security headers. A fake stands in for Nominatim, so the tests never touch the internet.

## The API

```bash
# Reports in progress, newest first (descriptions are never included)
curl https://localhost:7115/api/reports?status=inProgress

# One report and its public history
curl https://localhost:7115/api/reports/SL-7K4M2Q

# Every report with a pin, as GeoJSON for Leaflet, QGIS or an open data portal
curl https://localhost:7115/api/reports.geojson

# Report a fault, with an optional map pin
curl -X POST https://localhost:7115/api/reports \
  -H "Content-Type: application/json" \
  -d '{"streetName":"Garratt Lane","landmark":"Opposite the bus garage","faultType":"lightOut","latitude":51.4522,"longitude":-0.1948}'
```

There are more examples on the app's `/developers` page and in
[`StreetlightReports.http`](src/StreetlightReports/StreetlightReports.http). The OpenAPI document is at `/openapi/v1.json`.

## Project structure

```text
src/StreetlightReports/
├── Program.cs            Services, middleware and endpoints: the whole app wiring on one page
├── Domain/               FaultReport, StatusChange, MapPin, the service area and the status rules
├── Data/                 AppDbContext, migrations and the demo data seeder
├── Services/             The input model (validation rules), FaultReportService, queries and the Nominatim street finder
├── Api/                  Minimal API endpoints, the JSON shapes and GeoJSON
├── Pages/                Razor Pages: the resident journey, the staff area (queue, map, report) and error pages
├── Infrastructure/       Security headers, rate limiting, map settings, error pages, dates and form helpers
├── PixelArt/             The sprite library and the <pixel-sprite> tag helper
└── wwwroot/              CSS, JavaScript (site.js, maps.js), Leaflet, fonts and the favicon
tests/StreetlightReports.Tests/
docs/                     Learning guide and screenshots
```

## Roadmap

Built in small iterations:

1. ~~**Iteration 1:** report form, confirmation, staff queue with sign-in, JSON API.~~ Done.
2. ~~**Iteration 2: maps.** Pins and "use my location" on the form, a staff map, mini maps,
   a suggested street name, an "already reported" check and a GeoJSON layer.~~ Done.
3. **Photo uploads.** Optional photo with type and size checks, location metadata stripped,
   and files stored outside `wwwroot`.
4. **Email updates.** An optional email address for "fixed" notifications, with clear consent
   and a retention period.
5. **Partner API.** Authenticated endpoints (API keys or OAuth) so a lighting contractor's
   system can update statuses, with versioning.
6. **Also considered:** a "check the status of a report" page, real borough boundaries instead of
   a rectangle (SQL Server's geography type or PostGIS), SQL Server with an Azure deployment,
   and GitHub Actions CI.

## Learning notes

[`docs/learning-guide.md`](docs/learning-guide.md) explains how the app works step by step,
comparing each part with its Laravel equivalent and including the SQL that EF Core generates.
Section 18 covers the maps iteration.

## Author

Made by Ryan Lucas ([rlucas2100](https://github.com/rlucas2100)).
