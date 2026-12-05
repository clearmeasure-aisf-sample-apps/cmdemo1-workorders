# Exception tracking

What is guaranteed, and how `ExceptionTrackingTests` proves it.

## Guarantee

An unhandled exception on a machine-client (API) path returns **500** with `problem+json`:

- `type`, `status` (`500`), and a `traceId` are present in the body.
- The exception's **message** and **stack** are **not** leaked outside `Development` (the body contains neither the secret message nor any `at ...` stack frame).
- The exception is recorded **exactly once** by `Microsoft.AspNetCore.Diagnostics.ExceptionHandlerMiddleware`: one `aspnetcore.diagnostics.exceptions` measurement tagged `error.type=System.InvalidOperationException`. The same middleware writes one `Error` log, which the Azure Monitor distro exports as one `exceptions` row (with production log levels; `appsettings.json` keeps `Microsoft.AspNetCore` at `Warning`).

ASP.NET Core's problem-details writer already adds `traceId`; no production change is required.

## How `ExceptionTrackingTests` proves it

`src/IntegrationTests/Api/ExceptionTrackingTests.cs` builds the UI server with a throwing `IBus` and a capturing `ILoggerFactory`:

- `GET /api/diagnostics` returns **500**; the body parses as JSON with non-empty `type`, `status == 500`, and non-empty `traceId`.
- The body does **not** contain the secret message (`boom-secret`) and does **not** contain any `   at ` stack frame.
- Exactly **one** `aspnetcore.diagnostics.exceptions` measurement with `error.type` `System.InvalidOperationException` is recorded (a `MeterListener` on the `Microsoft.AspNetCore.Diagnostics` meter). The test asserts the metric, not the log, because `appsettings.Testing.json` lowers `Microsoft.AspNetCore` logging to `Critical`. A manual run with a capturing `ILoggerFactory` showed exactly one `Error` log from `ExceptionHandlerMiddleware` for the request.

## From traceId to the exceptions row

The body's `traceId` is a W3C id of the form `00-<traceid>-<spanid>-01`; `operation_Id` is the middle (`<traceid>`) part. To pull the matching row:

```kql
exceptions | where operation_Id == "<trace id part of traceId>"
```

## The two KQL files

- `scripts/appinsights/exceptions-new-types.kql` — exception types (`type`, `problemId`, `outerMessage` truncated to 120 chars) seen in the last 24h that were not seen in the 7 days before, with count and first seen.
- `scripts/appinsights/exceptions-by-operation.kql` — top 20 `problemId` by count over 24h, joined to `requests` on `operation_Id` to show the request name.

## Bugs found

None (verified against unmodified production code).

## Findings

- The in-process health check also logs an `Error` when its dependency throws, so one failing dependency can produce an `exceptions` row per health probe as well as per request. This is an observation, not a bug.
