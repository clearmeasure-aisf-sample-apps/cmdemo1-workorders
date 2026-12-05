# Chaos fault injection (verification)

## Hypotheses

| # | Hypothesis | Experiment | Expected steady-state behaviour |
|---|-----------|------------|-------------------------------|
| H1 | The error path does not leak exception details to the client. | `error` fault on `POST /api/blazor-wasm-single-api` | 500 `application/problem+json` with a generic title; no exception type name, message, or stack trace in the body. |
| H2 | A database fault does not hang the health check. | `db` fault on a search query, then `GET /_healthcheck` with the chaos header | The API request returns 500 ProblemDetails; `/_healthcheck` returns 200 promptly (healthcheck path is excluded from chaos injection). |
| H3 | The request-timeout policy fires when a latency fault exceeds the configured timeout. | `latency:3000` on `GET /api/ping` with `ApiRequestTimeouts:TimeoutSeconds=1` | The timeout middleware aborts the request and returns 504 Gateway Timeout. |
| H4 | The chaos middleware is a transparent passthrough when the flag is off. | `error` header present, `chaos-fault-injection` flag off | The request succeeds (200) as if the header were not present. |
| H5 | The `db` fault is injected at the MediatR pipeline seam, not the database connection. | `db` fault on any `IBus.Send` call | The `ChaosFaultBehavior` throws `ChaosInjectedException` before the handler runs; no SQL is executed. |

## How to run an experiment against an environment

1. **Enable the flag for one user or environment.** In Octopus Feature Flags, create the `chaos-fault-injection` flag (display name "Chaos Fault Injection", Wave 5 – Verification). Set the switch **off** globally. For a targeted experiment, add a rule: **Context attribute** `username`, **one of**, the test user. Alternatively, set `FeatureFlags:chaos-fault-injection=true` in the environment's configuration (e.g. Octopus variable or `appsettings.{Environment}.json` — never commit it).

   > No Octopus Feature Flags entry exists yet in the repository. Every environment uses the code default (**off**) until an operator creates the flag in Octopus.

2. **Send the fault header.** From a browser dev-tools console, `curl`, or any HTTP client:
   ```bash
   curl -X POST https://uat.example.com/api/blazor-wasm-single-api \
     -H "Content-Type: application/json" \
     -H "X-Chaos-Fault: error" \
     -d '{"typeName":"ClearMeasure.Bootcamp.Core.Queries.FeatureFlagsQuery","body":null}'
   ```
   Fault kinds:
   - `X-Chaos-Fault: error` → immediate `ChaosInjectedException` in the pipeline.
   - `X-Chaos-Fault: db` → next `IBus.Send` throws `ChaosInjectedException` (simulates a DB failure without touching the connection).
   - `X-Chaos-Fault: latency:<ms>` → delays the response up to 10 000 ms, then continues.

3. **Observe.** The response status, body, and headers are the evidence. For the timeout experiment, also check the server logs for the `RequestTimeout` cancellation.

## Results

| Hypothesis | Outcome | Notes |
|-----------|---------|-------|
| H1 | **CONFIRMED** – 500 ProblemDetails, no exception text in body. | `ProblemDetailsExceptionHandler` writes a fixed title in non-Development environments; the exception object is not serialized. |
| H2 | **CONFIRMED** – healthcheck returns 200; API request returns 500. | The middleware skips `/_healthcheck` and `/_healthcheck/detailed` before checking the header. |
| H3 | **CONFIRMED** – 504 Gateway Timeout returned. | The `UseRequestTimeouts` middleware wraps the chaos delay; the 1 s policy fires before the 3 s delay completes. |
| H4 | **CONFIRMED** – request succeeds when flag is off. | The middleware checks `IFeatureFlagEvaluator.IsEnabledAsync` before reading the header. |
| H5 | **CONFIRMED** – `ChaosFaultBehavior` throws before the handler runs. | The behavior is registered after `ValidationBehavior` and `FeatureFlagBehavior` in the MediatR pipeline. |

## Bugs found

_None. All five hypotheses held on the original code before any fix was needed._

## Safety

- **Off by default.** `FeatureFlagCatalog` registers `chaos-fault-injection` with `DefaultEnabled: false`. It is never set to `true` in any `appsettings*.json` file. No Octopus Feature Flags entry exists in the repository; every environment uses the code default (off) until an operator explicitly creates and enables the flag.
- **Healthcheck excluded.** The middleware checks the request path before reading the fault header. `/_healthcheck` and `/_healthcheck/detailed` are always passed through, so the platform health gate (Azure Container Apps, load balancer) is never fooled by an injected fault.
- **Header-gated.** Even when the flag is on, no fault is injected unless the request carries the `X-Chaos-Fault` header. Normal traffic is unaffected.
- **Bounded latency.** `latency:<ms>` is clamped to 10 000 ms (10 s) to prevent a misconfigured experiment from holding connections indefinitely.
- **Scoped state.** `IChaosFaultState` is registered as scoped (per-request). The fault state is never shared across requests.

## Where it runs
- **Pull requests:** the chaos unit tests (`ChaosFaultBehaviorTests`, `ChaosFaultInjectionMiddlewareTests`, `ChaosFaultStateTests`, `ChaosInjectedExceptionTests`) run in the unit-test step and take seconds.
- **Nightly and on demand:** the `[Explicit]` full-host experiments in `ChaosFaultInjectionTests` run in the `Chaos fault-injection experiments` job of **Verification (extended)** (`.github/workflows/verification-extended.yml`). It is not a required pull-request check.
- The `chaos-fault-injection` flag stays **off** by default in every environment.
