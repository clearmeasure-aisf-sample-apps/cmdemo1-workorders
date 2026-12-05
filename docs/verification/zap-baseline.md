# OWASP ZAP baseline scan (DAST)

An unauthenticated spider plus PASSIVE scan only (no active attacks), run against a LOCALLY started app.
`scripts/zap/Invoke-ZapBaseline.ps1` refuses any target other than 127.0.0.1/localhost/::1. Never point it at a
deployed environment.

## Prerequisites

- Java 17+ and the cross-platform ZAP package (tested with ZAP 2.17.1 + JDK 21).
- Release build of the solution.

## How to run

```powershell
dotnet build src/ChurchBulletin.sln -c Release
ZAP_HOME=<zap dir> pwsh scripts/zap/Invoke-ZapBaseline.ps1 -JavaHome <jdk dir> [-FailOn High|Medium|Low]
```

The script starts UI.Server on http://127.0.0.1:5090 (Development, temp SQLite DB), runs the Automation Framework
plan `scripts/zap/zap-baseline-plan.yaml` (requestor for /api/ping and /_healthcheck, spider 2 min, passive-scan
wait, JSON + Markdown report), prints alerts by risk, stops the server, and exits 1 when any alert at or above
`-FailOn` (default High) is not listed in `scripts/zap/accepted-alerts.json` (array of `{ "pluginId": "...",
"reason": "..." }`). Reports are copied to `scripts/zap/results/` (gitignored).

Tip: set `LocalTelemetry__LogDirectory` to a temp dir so Development telemetry files do not land in bin.

## Results (local run, 2026-12-03)

Before the fix (master code), spider found 21 URLs:

| Risk | Plugin | Alert | Instances |
|---|---|---|---|
| Medium | 10038 | Content Security Policy (CSP) Header Not Set | 2 |
| Medium | 10020 | Missing Anti-clickjacking Header | 2 |
| Low | 10021 | X-Content-Type-Options Header Missing | 5 |
| Informational | 10109 | Modern Web Application | 2 |
| Informational | 10050 | Retrieved from Cache | 2 |

After the fix (this branch), with `-FailOn Medium`:

| Risk | Plugin | Alert | Instances |
|---|---|---|---|
| Medium | 10055 | CSP: Failure to Define Directive with No Fallback | 2 |
| Medium | 10055 | CSP: Wildcard Directive | 2 |
| Medium | 10055 | CSP: script-src unsafe-inline | 2 |
| Medium | 10055 | CSP: style-src unsafe-inline | 2 |
| Informational | 10109 | Modern Web Application | 2 |
| Informational | 10050 | Retrieved from Cache | 1 |

With the default `-FailOn High` the scan passes (no High alerts).

## Bugs found

Missing browser hardening headers (reproduced on master): no code path set X-Content-Type-Options, X-Frame-Options
or any frame-ancestors policy (only /api/ping set nosniff), so the HTML shell and static files could be
MIME-sniffed and framed (clickjacking). Fixed by `src/UI/Server/Middleware/SecurityHeadersMiddleware.cs` (nosniff,
X-Frame-Options DENY, Content-Security-Policy frame-ancestors 'none'), registered first in
UseTransportAndStaticFiles; unit tests in `src/UnitTests/UI.Server/Middleware/SecurityHeadersMiddlewareTests.cs`.
ZAP alerts 10020 and 10021 disappear after the fix.

## Findings (not fixed)

A full Content-Security-Policy (default-src, script-src, style-src) is still missing; ZAP 10055 now flags the
frame-ancestors-only policy. A full policy for Blazor WebAssembly needs 'wasm-unsafe-eval' and has to cover the
inline scripts in UI/Client/wwwroot/index.html and the chat/AI script, so it should be designed and tested on its
own. "Retrieved from Cache" is informational. The scan is unauthenticated, so signed-in pages are only covered by
their shell.

## Limits

Passive only, unauthenticated, spider follows links in HTML only (Blazor WASM renders links client-side, so few
routes are discovered; the dynamic-exploration crawler covers signed-in routes).
