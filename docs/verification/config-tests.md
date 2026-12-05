# Verification technique: config tests

## What the technique verifies

Two properties of configuration binding, both checked at **startup** (never deferred to a live request):

1. **Present and valid.** The shipped defaults for every bound options section validate cleanly, and every
   `appsettings*.json` section in the repo validates against the options type it binds to.
2. **Fail fast with a clear message.** An invalid setting (zero, negative, or otherwise out of range) makes the
   host **throw `OptionsValidationException` during startup**, and the exception message **names the offending
   property**. Without `ValidateOnStart`, an invalid value is accepted at startup and only blows up — or silently
   disables a protection — when a real request arrives.

## How it works

Each options class in `src/UI/Server` (and `src/LlmGateway`) is registered with:

```csharp
services.AddOptions<TOptions>()
    .Bind(config.GetSection(TOptions.SectionName))
    .ValidateDataAnnotations()   // [Range(...)] attributes on the properties
    .ValidateOnStart();          // runs validation during host startup
```

Numeric properties that are nonsensical at zero/negative carry `[Range(1, int.MaxValue)]` (or `long.MaxValue`).
Where zero is documented as meaningful (e.g. `ApiRateLimitingOptions.QueueLimit` — 0 means "fail immediately"),
the range is `[Range(0, int.MaxValue)]`. Defaults are unchanged.

Cross-field / non-attribute rules get a dedicated `IValidateOptions<T>` implementation:

- `src/UI/Server/AutoReformatOptionsValidator.cs` — `PollInterval` and `ErrorRetryDelay` must be > 0.
- `src/LlmGateway/LlmHealthCheckOptionsValidator.cs` — `CacheDuration` must be > 0.

## Which options are validated

| Options type | Section | Validated rules |
|---|---|---|
| `ApiRateLimitingOptions` | `ApiRateLimiting` | `PermitLimit` ≥ 1, `WindowSeconds` ≥ 1, `SegmentsPerWindow` ≥ 1, `QueueLimit` ≥ 0 (0 = fail immediately) |
| `LlmRequestThrottleOptions` | `LlmRequestThrottle` | `MaxPromptChars` ≥ 1, `MaxChatHistoryEntries` ≥ 1, `MaxChatHistoryChars` ≥ 1, `PermitLimit` ≥ 1, `WindowSeconds` ≥ 1 |
| `ApiRequestTimeoutOptions` | `ApiRequestTimeouts` | `TimeoutSeconds` ≥ 0 (0 = no timeout policy) |
| `RequestBodyBufferingOptions` | `RequestBodyBuffering` | `BufferThreshold` ≥ 1 |
| `RequestDecompressionBombGuardOptions` | `RequestDecompressionBombGuard` | `MaxDecompressedBytes` ≥ 1 |
| `CsvImportRowLimitOptions` | `CsvImportRowLimit` | `MaxRows` ≥ 1 |
| `IdempotencyOptions` | `Idempotency` | `CacheEntrySeconds` ≥ 1, `MaxKeyLength` ≥ 1 |
| `ApiKeyAuthenticationOptions` | (bound section) | validates at startup (no numeric range) |
| `ServerCorsOptions` | (bound section) | validates at startup (no numeric range) |
| `AutoReformatOptions` | `AutoReformat` | `PollInterval` > 0, `ErrorRetryDelay` > 0 (`AutoReformatOptionsValidator`) |
| `LlmHealthCheckOptions` | `LlmHealthCheck` | `CacheDuration` > 0 (`LlmHealthCheckOptionsValidator`) |

## Tests

All in `src/UnitTests/UI.Server/Configuration` (namespace `ClearMeasure.Bootcamp.UnitTests.UI.Server.Configuration`):

- **`OptionsValidationTests.cs`** — for each bound type, the shipped defaults start a bare host without throwing;
  a `[Test]` per invalid value (0 / negative) starts the host and asserts the `OptionsValidationException` message
  names the property.
- **`AppSettingsValidationTests.cs`** — loads `src/UI/Server/appsettings.json` and every sibling `appsettings.*.json`
  from the repo path and asserts each options section validates against its options type.
- **`StartupFailsOnInvalidConfigTests.cs`** — starts the server host with an invalid value (e.g.
  `ApiRateLimiting:PermitLimit=0`) via in-memory config and asserts startup throws `OptionsValidationException`.

## How to run

```
dotnet test src/UnitTests -c Release --filter "FullyQualifiedName~UI.Server.Configuration"
```

## Findings (hardening; no reproduced bug)

Checked against the original code (`origin/master`): starting the server with `ApiRateLimiting:PermitLimit=0` and
`WindowSeconds=0` succeeds and `GET /api/ping` still returns 200, because the original code **silently clamps** most
nonsensical values (`SlidingWindowRule` uses `Math.Max(1, ...)`; body buffering, the decompression guard, idempotency and
the CSV row cap clamp too; a request timeout of 0 means "no timeout"). So invalid settings did not crash, but they were
accepted without a word and replaced by a different value than the one configured. The values that were not clamped are
the auto-reformat delays (`AutoReformat:PollIntervalSeconds` / `ErrorRetryDelaySeconds`; 0 makes the background loop
poll the database without pausing) and `LlmHealthCheck:CacheDuration`.

**Change.** Added `[Range(...)]` data-annotation attributes to every nonsensical-at-zero/negative numeric property
(defaults unchanged) and switched the registrations to
`AddOptions<T>().Bind(section).ValidateDataAnnotations().ValidateOnStart()`. Cross-field rules use dedicated
`IValidateOptions<T>` implementations. Invalid config now fails at startup with a message naming the property.
