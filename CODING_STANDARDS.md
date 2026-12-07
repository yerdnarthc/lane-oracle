# Coding Standards

Judgement-call review rules for LaneOracle. Mechanical checks (formatting, compilation warnings, trim analysis, unit tests, and Playwright E2E) live in CI and `.husky/pre-commit` rather than here.

## C# JSON Input DTOs

- Use `required` or nullable properties on validated JSON input DTOs instead of default-constructed `new()` objects or zero-valued enums, so omitted JSON fields fail validation instead of silently passing with a default value.

## HTTP Clients & Retries

- In retry loops over `HttpClient`, treat `TaskCanceledException` when `!cancellationToken.IsCancellationRequested` as a transient request timeout: retry with backoff and wrap exhausted attempts in the client's domain exception.
- When caching conditional HTTP validators (`ETag`, `Last-Modified`), drop stale validators if a `200 OK` response returns changed bytes without fresh validator headers. When prior manifest metadata is absent, compare against the on-disk content hash before overwriting existing files.

## Blazor UI & CSS Motion

- Keep `animation-duration: 0.01ms !important` global under `@media (prefers-reduced-motion: reduce)` while scoping `120ms` non-spatial color/opacity transitions separately so every animation class stays reduced-motion safe.
- Keep sticky above-the-fold onboarding stages (`--lo-stage: 0` and `1`) at `--lo-enter-y: 0px` and never apply `backdrop-filter` over `#draft-shader-canvas`.
- Keep normal-sized text on `text-gb-muted` (`#a89984`) or brighter (`>= 4.5:1`), reserving `text-gb-dim` (`#928374`) for non-text accents.
