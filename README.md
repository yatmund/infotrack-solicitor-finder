# InfoTrack — Conveyancing Solicitor Finder

A small full-stack app that automates extracting conveyancing solicitor contact details by
location from [solicitors.com](https://www.solicitors.com/conveyancing.html), and turns the
results into a sales-oriented insight report.

Built as a **.NET Core Web API + React/TypeScript SPA**, orchestrated with **.NET Aspire**.

> This is an intentionally over-engineered take-home: the scraping itself is deliberately
> dependency-free (no HTML-parsing libraries), while everything around it — orchestration,
> persistence, telemetry, error handling, testing — is built to a production bar.

---

## What it does

1. You give it a list of locations (seeded with the 8 from the brief: London, Birmingham,
   Leeds, Manchester, Sheffield, Bradford, Liverpool, Bristol) and can edit the list in the UI.
2. For each location it requests the conveyancing results page and **parses the HTML by hand**
   to extract each firm's name, address, phone, rating, review count, accreditations, and website.
3. It **upserts** firms into PostgreSQL (one row per firm, keyed by location + name) and produces a
   **standardised report**: per-location breakdowns, national "top rated" and "most reviewed" league
   tables, accreditation coverage, and — via each firm's first-seen timestamp — **newly appearing
   solicitors** (fresh sales leads). No duplicate snapshots accumulate.
4. On startup, a **background service seeds the database automatically** by scraping **every city
   the directory advertises** (≈21 UK cities, discovered at runtime — not just the brief's 8), so
   the app has data the moment you open it (see below). The UI also has an **"Add all UK cities"**
   button to search the full set on demand. After the initial seed it keeps **monitoring on a
   schedule** (every 15 min by default) and **alerts** — in-app (🔔 live via Server-Sent Events)
   and optionally to a webhook (Slack/Discord) — whenever a newly-appearing solicitor is detected.
5. **Smart search** (optional, fully local): a natural-language search that ranks firms by *meaning*
   rather than keywords, using on-device embeddings + PostgreSQL `pgvector`. Open it from the
   ✨ icon in the header. See [Smart search](#smart-search-local-semantic-search) below.

### Scraping pipeline & startup seeding

Scraping runs through a `System.Threading.Channels` producer/consumer pipeline
([`ChannelLocationScraper`](src/InfoTrack.Core/Scraping/ChannelLocationScraper.cs)): locations are
written to a channel and drained by a **bounded pool of worker tasks**, so concurrent outbound
requests are capped no matter how many locations are requested, and a single failing location is
logged and skipped rather than failing the run.

A hosted [`DatabaseSeeder`](src/InfoTrack.Api/Hosting/DatabaseSeeder.cs) `BackgroundService` runs
this pipeline on startup. By default it seeds **every city the directory lists** —
[`ILocationCatalog`](src/InfoTrack.Core/Scraping/ILocationCatalog.cs) discovers them at runtime
from the site's key-locations page (falling back to the default list if discovery fails). It runs
off the request path (never blocks the host), is fault-tolerant, and **skips if data already
exists**, so restarts are cheap.

**Speed:** the HTTP client requests gzip/brotli and decompresses transparently (the results pages
are ~120 KB raw) and reuses pooled connections; the channel worker pool defaults to 8 concurrent
locations. Both are tunable via configuration.

### How the site is scraped

The search form POSTs to `/prepare-search.asp` and 302-redirects to a clean URL of the form
`conveyancing+{location}.html`. The app resolves that URL directly. Each firm is a
`<div class="result-item">` block; the parser locates blocks by balanced-tag matching and pulls
fields out with small, explicit, unit-tested string operations (see
[`SolicitorsComHtmlParser`](src/InfoTrack.Infrastructure/Scraping/SolicitorsComHtmlParser.cs)
and [`Html`](src/InfoTrack.Infrastructure/Scraping/Html/Html.cs)).

### Smart search (local semantic search)

An optional, **fully local / GPU-free** semantic search ranks stored firms by relevance to a
plain-English query (e.g. *"firm experienced with new-build leasehold"*). It needs **no API keys,
no cloud calls, and no LLM** — embeddings run on the CPU in-process:

- **Embeddings** — [`all-MiniLM-L6-v2`](https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2)
  (384-dim) via `Microsoft.ML.OnnxRuntime` + `Microsoft.ML.Tokenizers`
  ([`OnnxEmbeddingGenerator`](src/InfoTrack.Infrastructure/SemanticSearch/OnnxEmbeddingGenerator.cs)).
  The model + vocab are fetched **once** into a local cache (a few ms per query thereafter).
- **Vector store** — a `vector(384)` column on `solicitors` with an **HNSW** cosine index; queries
  use `ORDER BY embedding <=> :query` via `pgvector`
  ([`PgVectorSemanticSearch`](src/InfoTrack.Infrastructure/SemanticSearch/PgVectorSemanticSearch.cs)).
- **Document** — each firm is embedded from its directory fields only (`Name — Location.
  Description. Accreditations: …`); in keeping with the project's no-HTML-parsing-library rule,
  there is **no external-site crawling**.
- **Indexing** — when enabled, the startup seeder backfills embeddings for any rows that lack one
  ([`SemanticIndexer`](src/InfoTrack.Infrastructure/SemanticSearch/SemanticIndexer.cs)); the
  `POST /api/search/semantic/reindex` endpoint triggers the same pass on demand.
- **Graceful degradation** — if the model can't be loaded (or nothing is indexed yet),
  `POST /api/search/semantic` transparently falls back to a keyword (ILIKE) filter, so the endpoint
  always returns ranked matches. The UI labels which mode produced the results.
- **Structured filters** — embeddings rank by *meaning*, not numbers, so constraints like rating and
  location are applied as real SQL (`WHERE Stars <= 3`, `ILIKE location`) *alongside* the semantic
  ranking. The panel exposes a location box and a rating filter; the free-text box is for the topic
  (e.g. "good for first-time buyers"), not for numeric constraints (typing "3 stars and below" in it
  won't filter by rating — use the filter).

It's **on by default**; turn it off with the AppHost `enable-semantic-search` parameter (or
`SemanticSearch:Enabled=false`) — see [Configuration](#configuration). The first run downloads
~90 MB of model assets (once, cached thereafter); the integration-test host disables it.

---

## Tech stack

| Concern | Choice |
|---|---|
| Orchestration | .NET Aspire 13 (AppHost + ServiceDefaults, dashboard) |
| API | ASP.NET Core Minimal API (.NET 10) |
| Frontend | React 19 + TypeScript + Vite (`Aspire.Hosting.JavaScript` / `AddViteApp`) |
| Database | PostgreSQL 18 + `pgvector` (EF Core 10 + Npgsql, `text[]` arrays, `vector(384)` + HNSW) |
| Semantic search | Local CPU embeddings (`all-MiniLM-L6-v2` via ONNX Runtime + ML.Tokenizers), pgvector cosine ANN — no GPU, no API keys, no external scraping libs |
| Background work | `BackgroundService` + `System.Threading.Channels` bounded worker pool (scheduled `PeriodicTimer` re-scrape) |
| Notifications | New-solicitor alerts via Server-Sent Events (in-app 🔔) + optional outbound webhook (Slack/Discord/generic) |
| Telemetry | OpenTelemetry traces/metrics/logs → Aspire dashboard; custom spans (scrape/search/embed/index/notify); metrics also pushed to **Prometheus** + visualised in **Grafana** |
| Logging | High-performance source-generated `[LoggerMessage]` |
| Errors | `IExceptionHandler` → RFC 9457 ProblemDetails |
| Tests | TUnit + TestContainers (PostgreSQL 18) + `WebApplicationFactory` |
| Quality bar | Central Package Management, `TreatWarningsAsErrors`, .NET analyzers, NuGet security audit |

### Solution layout

```
src/
  InfoTrack.AppHost          Aspire orchestrator: Postgres 18 (pgvector) + API + Vite SPA +
                             Prometheus + Grafana (prometheus/ and grafana/ bind-mount config)
  InfoTrack.ServiceDefaults  Shared OpenTelemetry / health / resilience wiring
  InfoTrack.Api              Minimal API, exception handler, CORS, OpenAPI, DI composition
  InfoTrack.Core             Domain model, abstractions, pure ReportBuilder, search orchestrator,
                             semantic-search contracts (SemanticSearch/)
  InfoTrack.Infrastructure   Hand-written scraper + parser, EF Core persistence, local semantic
                             search (SemanticSearch/: ONNX embeddings, pgvector)
frontend/                    React + TypeScript SPA (Vite)
tests/
  InfoTrack.UnitTests        Parser (vs. real saved page), ReportBuilder, URL builder
  InfoTrack.IntegrationTests API + repository against a real PostgreSQL container
db/schema.sql                Reference DDL (the app also auto-creates the schema)
```

---

## Prerequisites

- [.NET SDK 10](https://dotnet.microsoft.com/download) (10.0.300+)
- [Node.js](https://nodejs.org/) 20+ (tested on 24) and npm
- [Docker Desktop](https://www.docker.com/products/docker-desktop/) **running** — Aspire uses it
  for the PostgreSQL 18 container, and the integration tests use TestContainers.

---

## Running it (recommended: one command via Aspire)

```bash
# once, to install SPA dependencies
cd frontend && npm install && cd ..

# start everything: Postgres 18 + API + SPA + dashboard
dotnet run --project src/InfoTrack.AppHost
```

The Aspire dashboard URL is printed in the console. From there you can open the **frontend**,
hit the **API**, and inspect **traces/logs/metrics** for each search. The database schema is
created automatically on first start (EF Core `EnsureCreated`) — **no manual DB setup needed**,
and the connection string is injected by Aspire (you don't configure it).

### Running without Aspire (API + SPA separately)

Start a PostgreSQL 18 instance and point the API at it. The connection string is read from the
configuration key **`ConnectionStrings:solicitors`** (e.g. environment variable
`ConnectionStrings__solicitors`):

```bash
docker run -d --name solicitors-db -e POSTGRES_PASSWORD=postgres -p 5432:5432 pgvector/pgvector:pg18

# API  (from repo root)
ConnectionStrings__solicitors="Host=localhost;Database=solicitors;Username=postgres;Password=postgres" \
  dotnet run --project src/InfoTrack.Api
# → note the http URL it prints, e.g. http://localhost:5080

# SPA  (in another terminal)
cd frontend
VITE_API_PROXY="http://localhost:5080" npm run dev
```

On Windows PowerShell, set the variables with `$env:ConnectionStrings__solicitors="…"` before the
`dotnet run`, and `$env:VITE_API_PROXY="…"` before `npm run dev`.

The SPA calls `VITE_API_URL` when set (Aspire), otherwise it uses a relative `/api` path that
Vite proxies to `VITE_API_PROXY` (default `http://localhost:5080`). CORS is open in Development.

---

## Tests

TUnit runs on the Microsoft.Testing.Platform, so run the test projects directly:

```bash
# Unit tests (fast, no Docker) — parser validated against the real saved London page
dotnet run --project tests/InfoTrack.UnitTests

# Integration tests (require Docker) — spins up PostgreSQL 18 via TestContainers
dotnet run --project tests/InfoTrack.IntegrationTests
```

---

## Configuration

`src/InfoTrack.Api/appsettings.json`:

- `SolicitorsCom:BaseAddress` / `SolicitorsCom:AreaOfLaw` — the source site and area-of-law slug.
- `Cors:AllowedOrigins` — array of allowed SPA origins (empty ⇒ any origin allowed, for dev).
- `ConnectionStrings:solicitors` — PostgreSQL connection (injected by Aspire when orchestrated).
- `Scraping:MaxDegreeOfParallelism` — max locations scraped concurrently (default 8).
- `Seeding:Enabled` / `Seeding:SkipIfDataExists` — control the seeding background service. `SkipIfDataExists`
  only affects the *initial* startup scrape; recurring cycles always scrape so new firms are detected.
- `Seeding:Scope` — `AllCities` (default; discovers every city from the directory) or `DefaultLocations`.
- `Seeding:Interval` — how often to re-scrape and check for new solicitors (default `00:15:00`).
  Set to `00:00:00` to run once on startup only.

### New-solicitor alerts (`Notifications`)

When a monitoring cycle upserts a firm that wasn't stored before, it raises an alert on every
configured channel:

- **In-app (always on):** the SPA's 🔔 subscribes to `GET /api/notifications/stream` (Server-Sent
  Events) and shows a toast + badge; `GET /api/notifications` returns recent history on load.
- **Webhook (optional):** set `Notifications:Webhook:Url` to a Slack / Discord / generic incoming
  webhook. The POST body carries both `text` (Slack) and `content` (Discord) plus the structured
  `newSolicitors` list. Empty ⇒ disabled. (Real SMTP email isn't wired yet — easy to add behind the
  same `INewSolicitorNotifier` if you want it.)

### Smart search (`SemanticSearch`)

- `SemanticSearch:Enabled` — master switch (**on by default**). When on, the startup seeder backfills
  embeddings and the ✨ search uses vector ranking; when off, `/api/search/semantic` still works but
  returns keyword matches. Under Aspire this is driven by the **`enable-semantic-search` parameter**
  (default `true` in the AppHost `appsettings.json`) — override with
  `Parameters__enable-semantic-search=false` or `--Parameters:enable-semantic-search false`.
- `SemanticSearch:IndexOnStartup` — backfill embeddings after seeding (default `true`).
- `SemanticSearch:DefaultLimit` / `MaxLimit` — result-count default / cap.
- `SemanticSearch:IndexingBatchSize` — rows embedded per batch during indexing.
- `SemanticSearch:Embedding:AllowDownload` — fetch the model/vocab if missing (default `true`). Set
  `ModelPath` / `VocabPath` to use local files, or `CacheDirectory` to change where they're cached.

## Observability

Everything emits OpenTelemetry traces, metrics, and logs, correlated by trace id:

- **Aspire dashboard** (URL printed on startup) — live traces/metrics/logs. Within a request,
  ASP.NET Core → EF/Npgsql → outbound HTTP → custom spans
  (`semantic-search`, `embed`, `semantic-index`, `notify`, `scrape-location`, `monitor-cycle`)
  all share one trace id; logs carry it too.
- **Prometheus** (`prom/prometheus`) — scrapes the API's Prometheus exporter at `/metrics` (fixed
  host port `9464`, via `host.docker.internal`) for persistent history beyond the dashboard. This is
  a separate exporter from the dashboard's OTLP, so it doesn't clash with `UseOtlpExporter`.
- **Grafana** (`grafana/grafana`) — anonymous-admin, with the Prometheus datasource pre-provisioned
  (`grafana/config/provisioning`). Open it from the dashboard's resource list; add panels in Explore
  or drop dashboard JSON into `src/InfoTrack.AppHost/grafana/dashboards`.

The Prometheus/Grafana containers only run under the AppHost; a standalone API run still exposes
`/metrics` and traces to any `OTEL_EXPORTER_OTLP_ENDPOINT` you configure.

## Database

The schema is created automatically at startup. A reference DDL script is in
[`db/schema.sql`](db/schema.sql) for manual provisioning. No seed data is required.

The database image is `pgvector/pgvector:pg18` (PostgreSQL 18 with the `pgvector` extension) so the
`vector(384)` embedding column and its HNSW index can be created. If you're reusing an **existing
data volume** from before this change, drop it so `EnsureCreated` can rebuild the schema with the
new column (`docker volume rm` the Aspire Postgres volume, or delete the persistent volume).

## Notes & trade-offs

- **No third-party HTML parser** — by design, to show the extraction logic. Everything else uses
  appropriate libraries.
- **Per-location resilience**: one failing location is logged and skipped; the rest still return.
- EF Core uses `EnsureCreated()` to keep "clone and run" friction-free. To evolve the schema with
  proper migrations, install `dotnet-ef` and switch the startup call to `Database.MigrateAsync()`
  (a design-time factory is already provided).
