# Real-user monitoring (RUM)

## What it is

Real-user monitoring records how the *actual* browser of *actual* visitors experiences the app:
time to first byte, DOM ready, window load, largest contentful paint and layout shift. Synthetic
checks (health endpoints, acceptance tests) measure the system from the server side or from a
scripted browser; RUM measures the numbers the user really sees, including network conditions,
device speed and browser rendering.

## What is collected

Per page load, one beacon with:

- `Route` — `location.pathname` only. **No query string, no user id, no cookies.**
- `TtfbMs` — time to first byte (navigation entry `responseStart`).
- `DomContentLoadedMs` — DOM content loaded (`domContentLoadedEventEnd`).
- `LoadMs` — window load event (`loadEventEnd`).
- `LcpMs` — largest contentful paint, last observed value.
- `Cls` — cumulative layout shift, sum of shifts without recent user input.

Any metric the browser could not measure is sent as `null`.

## How it works

1. `src/UI/Client/wwwroot/js/rum.js` (loaded from `index.html`) waits for `window load` plus 3
   seconds, then reads the performance entries and posts the beacon.
2. The beacon is sent with `navigator.sendBeacon('/_rum', ...)` — no fetch/XHR is used. While the
   flag is off the endpoint drops the beacon with 204 (not 404), so browsers log no console error
   and the acceptance crawler stays clean.
3. `POST /_rum` is only recorded while the feature flag `rum-beacon` is enabled; it is **off by
   default**. The server records OpenTelemetry histograms `rum.ttfb`, `rum.dom_content_loaded`,
   `rum.load`, `rum.lcp` and `rum.cls`, tagged with a *normalized* route (numeric ids replaced by
   `{id}`), so routes aggregate instead of fragmenting.

## Turning it on

Set the feature flag `FeatureFlags:rum-beacon=true` (see `docs/feature-flags.md`). No Octopus flag
entry exists yet; the flag is read from configuration on the server.

## Application Insights

p75 LCP per route:

```kusto
customMetrics
| where name == 'rum.lcp'
| summarize p75 = percentile(value, 75) by tostring(customDimensions.route)
```

The same query works for `rum.ttfb`, `rum.dom_content_loaded`, `rum.load` and `rum.cls`.

## Privacy

No user id, no query string, no cookies, no header values are sent. Only the pathname (normalized)
and five numeric timing/layout metrics. Nothing free-form or personal crosses the wire.

## Limits

- LCP and CLS require the PerformanceObserver API — Chromium only in practice; other browsers
  report `null` for those two metrics.
- No sampling is implemented; every page load sends one beacon (small JSON body).
- Metrics reflect the moment the page was loaded; background tabs and long-running pages are not
  continuously monitored (one sample per navigation, taken 3 seconds after load).
