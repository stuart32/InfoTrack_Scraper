# InfoTrack Solicitor Prospecting


## Prerequisites

- .NET 8 SDK
- Node.js 20+

## Running

From the repository root:

```bash
./run.sh
```

This restores packages, builds the solution, installs client dependencies, and starts both servers:

| | URL |
|---|---|
| SPA | http://localhost:5173 |
| API (Swagger) | http://localhost:5001/swagger |

Open the SPA, choose locations, and press **Scrape now**. No database or configuration is
required — scraped data is stored in a JSON file (`data/runs.json`) created on first run.

### With Docker

If you'd rather not install .NET/Node locally:

```bash
docker compose up --build
```

Same URLs; the data store lives inside the container.

### Tests

```bash
dotnet test
```

Parser tests run against saved HTML fixtures, so they're offline and deterministic.

## What it does

For a set of UK cities it fetches conveyancing-solicitor listings from two directories
(solicitors.com and thesolicitordirectory.co.uk), merges the same firm across both sources,
scores each firm as a sales lead, flags firms newly seen since the previous run, and presents
them in a sortable, filterable table with summary charts.

## How it works

The backend is a small layered solution:

- **Core** — domain models (`Firm`, `Branch`, `ParsedListing`…), interfaces, and pure helpers
  (name/postcode normalisation, content hashing, lead scoring).
- **Infrastructure** — site adapters, HTML parsing, the repositories, and derivation services.
- **Api** — controllers, response DTOs, and configuration.

A scrape flows as:

1. **Fetch + parse** — one adapter per source (`ISiteAdapter`) fetches each city's page and parses
   the result. Adapters run concurrently with a per-host request cap.
2. **Store raw** — each run's listings are appended to a JSON file behind `IRunRepository`. The raw
   listings are the only thing persisted.
3. **Derive on read** — firms and branches are built from the stored runs on request: listings are
   unioned across runs, grouped into firms by **normalised name** and into branches by
   **name + postcode** (which is how the same firm is matched across the two sources), then scored
   and ranked.
4. **Serve** — the API returns the derived firms plus summary figures, with CORS enabled for the SPA.

Sources are configured in `appsettings.json` (`SiteConfigs`) — base URL, URL template, page count,
throttle, enabled flag — so a source can be tuned or turned off without code changes.

## Project structure

```
src/
  InfoTrack.Core            domain models, interfaces, helpers
  InfoTrack.Infrastructure  adapters, parsing, store, derivation
  InfoTrack.Api             controllers, DTOs, configuration
tests/
  InfoTrack.Tests           xUnit tests + HTML fixtures
client/                     React + Vite + TypeScript SPA
```

## Notes and trade-offs

- **No database.** Persistence is a JSON file behind `IRunRepository`, with an in-memory
  implementation used in tests. Adding a database is straightforward — it's just another
  `IRunRepository` implementation — but at this volume of data a file is comfortably manageable to
  start with.
- **Firms and branches are derived on read**, not stored — they're rebuilt from the raw runs on
  each request, so the view is never stale and there's nothing to keep in sync. If we wanted to
  keep them over time (e.g. to track a firm's history), they could be persisted just as easily by
  materialising the derived view after each run.
- **The lead score biases towards multi-branch firms.** It's `rating × log(1 + reviews) ×
  branchCount`, with branch count as the base multiplier — so a firm with several offices ranks
  above an equally-rated single-branch firm. That's deliberate: from a seller's point of view a
  larger firm means more fee earners and more potential InfoTrack users, so it's likely the
  higher-value target. Rating and reviews then refine the ordering.
- **Cross-source matching is heuristic** (normalised name + postcode); firms whose names differ
  beyond punctuation/suffixes, or whose postcodes differ, may not merge.
- **solicitors.com returns a rotating sample** of basic listings per request. Rather than
  brute-forcing the endpoint with repeated hits, the design choice is one polite fetch per run and
  to let a city's coverage build up over roughly 5–10 scrapes via the cumulative union across runs.
