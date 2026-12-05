# Rate limiting 429 spike

## Symptoms
- `429` responses with `Retry-After` and `X-RateLimit-Remaining: 0` on `/api/*` (including `/api/ping` and chat endpoints).
- `X-RateLimit-Limit` and `X-RateLimit-Reset` headers present on allowed responses.
- A burst of client traffic or a stuck client retry loop trips the sliding-window limit (100 requests per 60 s by default).

## Impact
- Legitimate clients are temporarily rejected; the app itself is healthy.

## Triage
1. `curl -s -D - https://<env-host>/api/ping` — confirm 429 with `Retry-After` and read `X-RateLimit-Remaining`.
2. `curl -s https://<env-host>/_telemetry` — check whether request volume (`requests` counts) is genuinely spiking from many sources or one client.
3. Check the `ApiRequestTimeouts` / rate-limit configuration for `<env>`: is the permit limit intentionally low for this environment, or was a client configured to retry without backoff?

## Fix
- One abusive/stuck client -> tell that client to honour `Retry-After` and back off; no server change needed.
- Genuinely low limit for a busy environment -> raise the sliding-window permit limit in the environment's configuration and redeploy.
- LLM chat 429s specifically -> the chat route has its own throttle (`LlmRequestThrottleOptions`); tune its window, not the general API limit.

## Escalate
If the limit is correct and traffic is normal but 429s persist, raise an issue per [../support.md](../support.md) with the environment and header values.

## Related
- [ops/feature-flags.md](../ops/feature-flags.md) — rate limit applies to `/api/features/flags` probes too.
- [health-endpoints.md](../health-endpoints.md) — `/api/ping` probe semantics.
- [environments.md](../environments.md) — environment names for configuration lookup.
